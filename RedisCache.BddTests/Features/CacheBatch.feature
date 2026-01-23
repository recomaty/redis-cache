Feature: Cache batch operations
  Scenario: Execute a batch of operations
    Given a Redis cache
    When I execute a batch that sets integer 7 under key "cache:batch:int" and complex value with id 2 and name "beta" and active false under key "cache:batch:complex" and adds items "item-1" and "item-2" to list "cache:batch:list"
    Then getting integer under key "cache:batch:int" returns 7
    And getting complex value under key "cache:batch:complex" returns id 2 name "beta" and active false
    And list "cache:batch:list" contains items "item-1" and "item-2"
